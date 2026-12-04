using System;
using System.Linq;
using DevBetterWeb.Core.Entities;
using DevBetterWeb.Core.Events;
using Xunit;

namespace DevBetterWeb.UnitTests.Core.Entities.MemberTests;

public class MemberUpdateAddress
{
  private string _initialAddress = "";
  private string _initialCity = "";
  private string _initialCountry = "";
  private string _initialPostalCode = "";
  private string _initialState = "";

  private Member GetMemberWithDefaultAddress()
  {
    _initialAddress = Guid.NewGuid().ToString();
    _initialCity = Guid.NewGuid().ToString();
    _initialCountry = Guid.NewGuid().ToString();
    _initialPostalCode = Guid.NewGuid().ToString();
    _initialState = Guid.NewGuid().ToString();

    var member = MemberHelpers.CreateWithDefaultConstructor();
    member.UpdateAddress(_initialAddress);
    member.UpdateShippingAddress(_initialAddress, _initialCity, _initialState, _initialPostalCode, _initialCountry);
    member.ClearDomainEvents();

    return member;
  }

  [Fact]
  public void SetsAddress()
  {
    string newAddress = Guid.NewGuid().ToString();
    string newCity = Guid.NewGuid().ToString();
    string newCountry = Guid.NewGuid().ToString();
    string newPostalCode = Guid.NewGuid().ToString();
    string newState = Guid.NewGuid().ToString();

		var member = GetMemberWithDefaultAddress();
		member.UpdateAddress(newAddress);
		member.UpdateShippingAddress(newAddress, newCity, newState, newPostalCode, newCountry);

		Assert.Equal(newAddress, member.Address);
  }

  [Fact]
  public void RecordsEventIfAddressChanges()
  {
    string newAddress = Guid.NewGuid().ToString();
    string newCity = Guid.NewGuid().ToString();
    string newCountry = Guid.NewGuid().ToString();
    string newPostalCode = Guid.NewGuid().ToString();
    string newState = Guid.NewGuid().ToString();

		var member = GetMemberWithDefaultAddress();
		member.UpdateAddress(newAddress);
		member.UpdateShippingAddress(newAddress, newCity, newState, newPostalCode, newCountry);
		var eventCreated = (MemberHomeAddressUpdatedEvent)member.DomainEvents.First();

    Assert.Same(member, eventCreated.Member);
    Assert.Equal("Address", eventCreated.UpdateDetails);
  }

  [Fact]
  public void RecordsNoEventIfAddressDoesNotChange()
  {
    var member = GetMemberWithDefaultAddress();
		member.UpdateAddress(_initialAddress);
		member.UpdateShippingAddress(_initialAddress, _initialCity, _initialState, _initialPostalCode, _initialCountry);

		Assert.Empty(member.DomainEvents);
  }

  [Fact]
  public void RecordsShippingAddressEventWithPreviousAddress()
  {
    var member = GetMemberWithDefaultAddress();
    member.UpdateShippingAddress(_initialAddress, "London", _initialState, _initialPostalCode, _initialCountry);
    var eventCreated = member.DomainEvents.OfType<MemberAddressUpdatedEvent>().Single();

    Assert.NotNull(eventCreated.OldAddress);
    Assert.Equal(_initialCity, eventCreated.OldAddress!.City);
    Assert.Equal("London", member.ShippingAddress!.City);
    Assert.NotEqual(eventCreated.OldAddress.ToCityStateCountryString(), member.ShippingAddress.ToCityStateCountryString());
  }

  [Fact]
  public void RecordsShippingAddressEventWithNoPreviousAddressGivenFirstAddress()
  {
    var member = MemberHelpers.CreateWithDefaultConstructor();
    member.UpdateShippingAddress("", "Kent", "", "", "United States of America");
    var eventCreated = member.DomainEvents.OfType<MemberAddressUpdatedEvent>().Single();

    Assert.Null(eventCreated.OldAddress);
  }

  [Fact]
  public void RecordsEventWithAppendedDetailsIfOtherThingsChanged()
  {
    string newDiscord = Guid.NewGuid().ToString();

    var member = GetMemberWithDefaultAddress();
    member.UpdateName("kylo", "ren");
    member.UpdateDiscord(newDiscord);
    var eventCreated = (MemberUpdatedEvent)member.DomainEvents.First();

    Assert.Same(member, eventCreated.Member);
    Assert.Equal("Name,Discord Username", eventCreated.UpdateDetails);
  }
}
